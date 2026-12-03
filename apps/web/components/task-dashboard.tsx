import { Box, Button, Divider, Paper, Stack, TextField, Typography } from '@mui/material';
import type { TaskItem } from '../lib/contracts';

interface TaskDashboardProps {
  tasks: TaskItem[];
  createTaskAction: (formData: FormData) => Promise<void>;
  completeTaskAction: (formData: FormData) => Promise<void>;
  updateTaskAction: (formData: FormData) => Promise<void>;
  deleteTaskAction: (formData: FormData) => Promise<void>;
}

export function TaskDashboard({
  tasks,
  createTaskAction,
  completeTaskAction,
  updateTaskAction,
  deleteTaskAction
}: TaskDashboardProps) {
  return (
    <Stack spacing={3}>
      <Paper sx={{ p: 3 }}>
        <Stack spacing={2} component="form" action={createTaskAction}>
          <Typography variant="h6">Create task</Typography>
          <TextField label="Title" name="title" required inputProps={{ 'data-testid': 'task-title-input' }} />
          <TextField
            label="Description"
            name="description"
            multiline
            minRows={3}
            inputProps={{ 'data-testid': 'task-description-input' }}
          />
          <Button type="submit" variant="contained" data-testid="create-task-button">
            Add task
          </Button>
        </Stack>
      </Paper>
      <Paper sx={{ p: 3 }}>
        <Stack spacing={2}>
          <Typography variant="h6">Tenant tasks</Typography>
          {tasks.length == 0 ? (
            <Typography color="text.secondary">No tasks yet for this tenant.</Typography>
          ) : (
            tasks.map(task => (
              <Stack key={task.id} spacing={1.5} data-testid={`task-${task.id}`}>
                <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" gap={2}>
                  <Stack spacing={0.5} minWidth={0}>
                    <Typography variant="subtitle1" sx={{ overflowWrap: 'anywhere' }}>{task.title}</Typography>
                    <Typography color="text.secondary" sx={{ overflowWrap: 'anywhere' }}>
                      {task.description || 'No description provided.'}
                    </Typography>
                  </Stack>
                  <Stack alignItems={{ xs: 'flex-start', sm: 'flex-end' }} spacing={1}>
                    <Typography variant="body2" color="text.secondary">
                      {task.status}
                    </Typography>
                    {task.status !== 'Completed' ? (
                      <Stack component="form" action={completeTaskAction}>
                        <input type="hidden" name="taskId" value={task.id} />
                        <Button type="submit" variant="outlined" data-testid={`complete-task-${task.id}`}>
                          Mark complete
                        </Button>
                      </Stack>
                    ) : null}
                  </Stack>
                </Stack>
                <Box component="details">
                  <Typography
                    component="summary"
                    color="primary"
                    sx={{
                      alignItems: 'center',
                      cursor: 'pointer',
                      display: 'inline-flex',
                      minHeight: 44,
                      width: 'fit-content'
                    }}
                    data-testid={`task-details-${task.id}`}>
                    View details and edit
                  </Typography>
                  <Stack spacing={2} sx={{ mt: 2, pl: { sm: 2 } }}>
                    <Typography variant="body2" color="text.secondary">
                      Task ID: {task.id}
                    </Typography>
                    <Typography variant="body2" color="text.secondary">
                      Created {new Date(task.createdAtUtc).toLocaleString()} · updated {new Date(task.updatedAtUtc).toLocaleString()}
                    </Typography>
                    <Stack component="form" action={updateTaskAction} spacing={2}>
                      <input type="hidden" name="taskId" value={task.id} />
                      <TextField label="Title" name="title" required defaultValue={task.title} />
                      <TextField
                        label="Description"
                        name="description"
                        multiline
                        minRows={3}
                        defaultValue={task.description ?? ''}
                      />
                      <Button type="submit" variant="outlined" data-testid={`update-task-${task.id}`}>
                        Save changes
                      </Button>
                    </Stack>
                    <Box component="details">
                      <Typography
                        component="summary"
                        color="error"
                        sx={{
                          alignItems: 'center',
                          cursor: 'pointer',
                          display: 'inline-flex',
                          minHeight: 44,
                          width: 'fit-content'
                        }}>
                        Delete task
                      </Typography>
                      <Stack component="form" action={deleteTaskAction} spacing={1.5} sx={{ mt: 1.5 }}>
                        <input type="hidden" name="taskId" value={task.id} />
                        <Typography variant="body2" color="text.secondary">
                          This permanently removes the task for the current tenant.
                        </Typography>
                        <Button type="submit" color="error" variant="contained" data-testid={`delete-task-${task.id}`}>
                          Confirm delete
                        </Button>
                      </Stack>
                    </Box>
                  </Stack>
                </Box>
                <Divider />
              </Stack>
            ))
          )}
        </Stack>
      </Paper>
    </Stack>
  );
}
